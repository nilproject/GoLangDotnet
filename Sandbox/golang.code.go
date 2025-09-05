package main

import "fmt"
import "strconv"

func getStringWithNum() string {
	return "test" + strconv.Itoa(1);
}

func getStr(a int) string {
	if a == 1 {
		return "str1\n";
	} else {
		return "str2\n";
	}
}

func main() {
	fmt.Print(getStr(1))
	fmt.Print(getStr(2))
	fmt.Print(getStringWithNum())
}